using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Messaging.Commands
{
    [TestFixture]
    public class CommandQueueManagerFixture : CoreTest<CommandQueueManager>
    {
        [SetUp]
        public void Setup()
        {
            var id = 0;
            var commands = new List<CommandModel>();

            Mocker.GetMock<ICommandRepository>()
                  .Setup(s => s.Insert(It.IsAny<CommandModel>()))
                  .Returns<CommandModel>(c =>
                  {
                      c.Id = id + 1;
                      commands.Add(c);
                      id++;

                      return c;
                  });

            Mocker.GetMock<ICommandRepository>()
                  .Setup(s => s.Get(It.IsAny<int>()))
                  .Returns<int>(c =>
                  {
                      return commands.SingleOrDefault(e => e.Id == c);
                  });
        }

        [Test]
        public void should_not_remove_commands_for_five_minutes_after_they_end()
        {
            var command = Subject.Push<RefreshMonitoredDownloadsCommand>(new RefreshMonitoredDownloadsCommand());

            // Start the command to mimic CommandQueue's behaviour
            command.StartedAt = DateTime.Now;
            command.Status = CommandStatus.Started;

            Subject.Start(command);
            Subject.Complete(command, "All done");
            Subject.CleanCommands();

            Subject.Get(command.Id).Should().NotBeNull();

            Mocker.GetMock<ICommandRepository>()
                  .Verify(v => v.Get(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_queue_an_identical_command_only_once_within_one_batch()
        {
            var result = Subject.PushMany(new List<AuthorSearchCommand>
            {
                new AuthorSearchCommand { AuthorId = 7 },
                new AuthorSearchCommand { AuthorId = 7 }
            });

            result.Should().HaveCount(1);
            Mocker.GetMock<ICommandRepository>()
                  .Verify(v => v.InsertMany(It.Is<IList<CommandModel>>(c => c.Count == 1)), Times.Once());
        }

        [Test]
        public void should_queue_each_distinct_command_in_a_batch()
        {
            var result = Subject.PushMany(new List<AuthorSearchCommand>
            {
                new AuthorSearchCommand { AuthorId = 7 },
                new AuthorSearchCommand { AuthorId = 8 },
                new AuthorSearchCommand { AuthorId = 7 }
            });

            result.Select(c => ((AuthorSearchCommand)c.Body).AuthorId).Should().BeEquivalentTo(new[] { 7, 8 });
        }

        [Test]
        public void should_skip_a_command_that_is_already_queued()
        {
            Subject.PushMany(new List<AuthorSearchCommand> { new AuthorSearchCommand { AuthorId = 7 } });

            var result = Subject.PushMany(new List<AuthorSearchCommand> { new AuthorSearchCommand { AuthorId = 7 } });

            result.Should().BeEmpty();
        }
    }
}
